import { ValidationMessage } from 'Components/Form/FormInput';
import translate from 'Utilities/String/translate';
import { NamingExamples, NamingSettingsModel } from './useNamingSettings';

export type NamingFormat = keyof Pick<
  NamingSettingsModel,
  | 'hierarchicalChapterFormat'
  | 'chronologicalChapterFormat'
  | 'sequentialChapterFormat'
  | 'seriesFolderFormat'
  | 'editionFolderFormat'
  | 'volumeFolderFormat'
  | 'specialsFolderFormat'
>;

interface NamingFormatTexts {
  helpTexts: string[];
  errors: ValidationMessage[];
}

function addExample(
  texts: NamingFormatTexts,
  example: string | null,
  label: string,
  invalidMessage: string
) {
  if (example) {
    texts.helpTexts.push(`${label}: ${example}`);
  } else {
    texts.errors.push({ message: invalidMessage });
  }
}

function getNamingFormatTexts(
  examples: NamingExamples | undefined
): Record<NamingFormat, NamingFormatTexts> {
  const create = (): NamingFormatTexts => ({ helpTexts: [], errors: [] });
  const texts: Record<NamingFormat, NamingFormatTexts> = {
    hierarchicalChapterFormat: create(),
    chronologicalChapterFormat: create(),
    sequentialChapterFormat: create(),
    seriesFolderFormat: create(),
    editionFolderFormat: create(),
    volumeFolderFormat: create(),
    specialsFolderFormat: create(),
  };

  if (!examples) {
    return texts;
  }

  const singleChapter = translate('SingleChapter');
  const singleChapterInvalid = translate('SingleChapterInvalidFormat');
  const multiChapter = translate('MultiChapter');
  const multiChapterInvalid = translate('MultiChapterInvalidFormat');
  const example = translate('Example');
  const invalid = translate('InvalidFormat');

  addExample(
    texts.hierarchicalChapterFormat,
    examples.hierarchicalChapterExample,
    singleChapter,
    singleChapterInvalid
  );
  addExample(
    texts.hierarchicalChapterFormat,
    examples.multiChapterExample,
    multiChapter,
    multiChapterInvalid
  );
  addExample(
    texts.chronologicalChapterFormat,
    examples.chronologicalChapterExample,
    example,
    invalid
  );
  addExample(
    texts.sequentialChapterFormat,
    examples.sequentialChapterExample,
    singleChapter,
    singleChapterInvalid
  );
  addExample(
    texts.sequentialChapterFormat,
    examples.sequentialMultiChapterExample,
    multiChapter,
    multiChapterInvalid
  );
  addExample(
    texts.seriesFolderFormat,
    examples.seriesFolderExample,
    example,
    invalid
  );
  addExample(
    texts.editionFolderFormat,
    examples.editionFolderExample,
    example,
    invalid
  );
  addExample(
    texts.volumeFolderFormat,
    examples.volumeFolderExample,
    example,
    invalid
  );
  addExample(
    texts.specialsFolderFormat,
    examples.specialsFolderExample,
    example,
    invalid
  );

  return texts;
}

export default getNamingFormatTexts;
